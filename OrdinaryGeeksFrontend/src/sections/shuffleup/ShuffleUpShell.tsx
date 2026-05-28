import { Route, Routes } from 'react-router-dom';
import { GamePickerPage } from './pages/GamePickerPage';
import { LobbyPage } from './pages/LobbyPage';
import { TablePage } from './pages/TablePage';
import { SpadesLobbyPage } from './pages/SpadesLobbyPage';
import { SpadesTablePage } from './pages/SpadesTablePage';
import { HeartsLobbyPage } from './pages/HeartsLobbyPage';
import { HeartsTablePage } from './pages/HeartsTablePage';
import { GinRummyLobbyPage } from './pages/GinRummyLobbyPage';
import { GinRummyTablePage } from './pages/GinRummyTablePage';
import { PokerLobbyPage } from './pages/PokerLobbyPage';
import { PokerTablePage } from './pages/PokerTablePage';
import './shuffleup.css';

export function ShuffleUpShell() {
  return (
    <Routes>
      <Route index element={<GamePickerPage />} />
      <Route path="blackjack" element={<LobbyPage />} />
      <Route path="blackjack/table/:tableId" element={<TablePage />} />
      <Route path="spades" element={<SpadesLobbyPage />} />
      <Route path="spades/table/:tableId" element={<SpadesTablePage />} />
      <Route path="hearts" element={<HeartsLobbyPage />} />
      <Route path="hearts/table/:tableId" element={<HeartsTablePage />} />
      <Route path="ginrummy" element={<GinRummyLobbyPage />} />
      <Route path="ginrummy/table/:tableId" element={<GinRummyTablePage />} />
      <Route path="poker" element={<PokerLobbyPage />} />
      <Route path="poker/table/:tableId" element={<PokerTablePage />} />
    </Routes>
  );
}
