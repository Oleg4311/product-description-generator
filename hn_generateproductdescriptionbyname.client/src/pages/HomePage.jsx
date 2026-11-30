import { useState, useEffect } from "react";
import { useDispatch, useSelector } from "react-redux";
import {
  Alert,
  AppBar,
  Toolbar,
  Box,
  Input,
  FormControl,
  Typography,
  Button,
  Paper,
  Table,
  TableBody,
  TableCell,
  TableRow,
  useMediaQuery,
  useTheme,
} from "@mui/material";
import { validateNotEmptyAndLength } from "../utils/validator";
import { fetchDataAsync, fetchStatusAsync } from "../features/dataSlice";
import CategoryModal from "../components/ui/Modal.jsx";

function HomePage() {
  const [inputValue, setInputValue] = useState("");
  const [errorMessage, setErrorMessage] = useState("");
  const [isModalOpen, setIsModalOpen] = useState(false);
  const dispatch = useDispatch();
  const theme = useTheme();
  const isMobile = useMediaQuery(theme.breakpoints.down("sm"));

  // Используем useSelector, чтобы получить статус загрузки и данные из Redux store
  const {
    status,
    result,
    error: fetchError,
    mode,
    categories,
    statusError,
  } = useSelector((state) => state.data);

  useEffect(() => {
    dispatch(fetchStatusAsync());
  }, [dispatch]);

  const handleInputChange = (event) => {
    const input = event.target.value;
    setInputValue(input);
    setErrorMessage(validateNotEmptyAndLength(input).message);
  };

  const search = async (query, category) => {
    const action = await dispatch(fetchDataAsync({ query, category }));
    // Категорию определить не удалось - сразу предлагаем выбрать вручную
    if (fetchDataAsync.fulfilled.match(action) && !action.payload.category) {
      setIsModalOpen(true);
    }
  };

  const handleSubmit = (event) => {
    event.preventDefault();
    const validationResult = validateNotEmptyAndLength(inputValue);
    if (!validationResult.isValid) {
      setErrorMessage(validationResult.message);
      return;
    }
    search(inputValue);
  };

  const handleApply = (category) => {
    setIsModalOpen(false);
    search(result.query, category);
  };

  const renderResult = () => {
    if (!result) {
      return null;
    }

    return (
      <Paper sx={{ p: 2, width: "100%", maxWidth: 600 }} data-testid="result">
        <Typography variant="h6" sx={{ overflowWrap: "anywhere" }}>{result.query}</Typography>
        {result.category && (
          <Typography sx={{ mb: 1 }}>Категория: {result.category}</Typography>
        )}
        {result.message && <Alert severity="info">{result.message}</Alert>}
        {result.characteristics.length > 0 && (
          <Table size="small">
            <TableBody>
              {result.characteristics.map((characteristic) => (
                <TableRow key={characteristic.name}>
                  <TableCell component="th" scope="row">{characteristic.name}</TableCell>
                  <TableCell>{characteristic.value}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        )}
        {result.sourceUrl && (
          <Typography variant="body2" sx={{ mt: 1, overflowWrap: "anywhere" }}>
            Источник: {result.mode === "stub" ? `${result.sourceUrl} (вымышленный адрес)` : result.sourceUrl}
          </Typography>
        )}
        <Button sx={{ mt: 1 }} onClick={() => setIsModalOpen(true)} disabled={categories.length === 0}>
          Выбрать другую категорию
        </Button>
      </Paper>
    );
  };

  return (
    <div>
      <AppBar>
        <Toolbar
          sx={{
            backgroundColor: "#2C2C2C",
          }}
        >
          <Typography
            variant="h6"
            component="h1"
            sx={{
              display: "flex",
              justifyContent: "center",
              textAlign: "center",
              flexGrow: 1,
              fontFamily: "Arial, sans-serif",
              color: "white", // Установите цвет, который лучше сочетается с фоном
            }}
          >
            Сервис генерации наименования и характеристик СТЕ в универсальном
            виде
          </Typography>
        </Toolbar>
      </AppBar>
      <Box
        sx={{
          display: "flex",
          flexDirection: "column",
          alignItems: "center",
          gap: 3,
          pt: 16,
          pb: 4,
        }}
      >
        {mode === "stub" && (
          <Alert severity="warning" variant="filled" sx={{ maxWidth: 600 }}>
            Демо-режим: внешние сервисы не подключены. Значения синтетические и не
            описывают введённый товар.
          </Alert>
        )}
        {statusError && <Alert severity="error">{statusError}</Alert>}
        <Box
          component="form"
          onSubmit={handleSubmit}
          sx={{
            display: "flex",
            flexDirection: isMobile ? "column" : "row",
            alignItems: "center",
            justifyContent: "center",
            gap: isMobile ? 2 : 0,
            width: "100%",
          }}
        >
          <FormControl variant="filled" sx={{ width: isMobile ? "100%" : 400 }}>
            <Input
              value={inputValue}
              onChange={handleInputChange}
              placeholder="Введите название товара"
              inputProps={{ "aria-label": "Название товара" }}
              sx={{ height: "56px", px: 1, bgcolor: "background.paper" }}
              error={Boolean(errorMessage)}
              fullWidth
            />
          </FormControl>
          <Button
            type="submit"
            variant="contained"
            color="primary"
            disabled={status === "loading"}
            sx={{
              height: "56px",
              width: isMobile ? "100%" : "auto",
              ml: isMobile ? 0 : "-1px",
            }}
          >
            Получить данные
          </Button>
        </Box>
        {errorMessage && <Alert severity="error">{errorMessage}</Alert>}
        {status === "loading" && <Typography>Загрузка...</Typography>}
        {status === "failed" && <Alert severity="error">{fetchError}</Alert>}
        {renderResult()}
        {isModalOpen && result && (
          <CategoryModal
            onClose={() => setIsModalOpen(false)}
            onApply={handleApply}
            mainCategory={result.categories[0]}
            closestCategories={result.categories.slice(1, 4)}
            allCategories={categories}
          />
        )}
      </Box>
    </div>
  );
}

export default HomePage;
