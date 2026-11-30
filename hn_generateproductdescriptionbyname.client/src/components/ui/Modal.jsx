import { useState } from 'react';
import { Box, Modal, Button, Checkbox, FormControlLabel, Select, MenuItem, Typography, MobileStepper, IconButton, Radio, RadioGroup } from '@mui/material';
import KeyboardArrowLeft from '@mui/icons-material/KeyboardArrowLeft';
import KeyboardArrowRight from '@mui/icons-material/KeyboardArrowRight';

// Выбор категории в три шага: определённая -> ближайшие -> все из справочника.
// Компонент монтируется заново при каждом открытии, поэтому состояние всегда чистое.
function CategoryModal({ onClose, onApply, mainCategory, closestCategories, allCategories }) {
    const [page, setPage] = useState(0);
    const [selected, setSelected] = useState('');

    const pages = [
        mainCategory && (
            <FormControlLabel
                key="main"
                control={<Checkbox checked={selected === mainCategory} onChange={(e) => setSelected(e.target.checked ? mainCategory : '')} />}
                label={mainCategory}
            />
        ),
        closestCategories.length > 0 && (
            <RadioGroup key="closest" value={selected} onChange={(e) => setSelected(e.target.value)}>
                {closestCategories.map(category => (
                    <FormControlLabel key={category} value={category} control={<Radio />} label={category} />
                ))}
            </RadioGroup>
        ),
        <Select key="all" fullWidth value={allCategories.includes(selected) ? selected : ''} onChange={(e) => setSelected(e.target.value)} displayEmpty inputProps={{ 'aria-label': 'Все категории' }}>
            <MenuItem value=""><em>Выберите опцию</em></MenuItem>
            {allCategories.map(category => (
                <MenuItem key={category} value={category}>{category}</MenuItem>
            ))}
        </Select>,
    ].filter(Boolean);

    const maxPages = pages.length;

    const goTo = (nextPage) => {
        setPage(nextPage);
        setSelected('');
    };

    return (
        <Modal open onClose={onClose}>
            <Box sx={{
                position: 'absolute', top: '50%', left: '50%', transform: 'translate(-50%, -50%)',
                bgcolor: 'background.paper', boxShadow: 24, p: 4,
                width: 'min(500px, 92vw)',
                maxHeight: '90vh', overflow: 'auto',
                display: 'flex', flexDirection: 'column',
            }}>
                <Typography variant="h6" sx={{ mb: 2 }}>Вы можете выбрать категорию и нажать Применить</Typography>
                {pages[page]}
                {maxPages > 1 && (
                    <>
                        <Typography variant="body1" sx={{ mt: 2 }}>Если среди предложенных вариантов нет вашей категории, продолжите выбор на другой странице</Typography>
                        <MobileStepper
                            variant="dots"
                            steps={maxPages}
                            position="static"
                            activeStep={page}
                            nextButton={
                                <IconButton size="small" aria-label="Следующая страница" onClick={() => goTo(page + 1)} disabled={page === maxPages - 1}>
                                    <KeyboardArrowRight />
                                </IconButton>
                            }
                            backButton={
                                <IconButton size="small" aria-label="Предыдущая страница" onClick={() => goTo(page - 1)} disabled={page === 0}>
                                    <KeyboardArrowLeft />
                                </IconButton>
                            }
                        />
                    </>
                )}
                <Button onClick={() => onApply(selected)} disabled={!selected} sx={{ mt: 2 }}>
                    Применить
                </Button>
            </Box>
        </Modal>
    );
}

export default CategoryModal;
